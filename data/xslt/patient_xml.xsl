<?xml version="1.0" encoding="UTF-8"?>
<xsl:stylesheet xmlns:xsl="http://www.w3.org/1999/XSL/Transform" xmlns:cb="http://www.univ-grenoble-alpes.fr/l3miage/medical" xmlns:act="http://www.univ-grenoble-alpes.fr/l3miage/actes" version="1.0" exclude-result-prefixes="cb act">
    <xsl:output method="xml"/>
    <!--  Pour la transformation XSLT qui génère la fiche XML d'un patient, on avait au départ deux versions qui
          tournaient bien et sortaient le même résultat : une première version jouait plus la carte des xsl:if pour tester 
          la présence de l'étage , du numéro de rue ou de l'intervenant , avec en plus l'indentation et l'encodage explicités sur xsl:output, 
          tandis qu'une seconde version découpait tout en petits templates ciblés (étage, numéro, @intervenant) déclenchés par xsl:apply-templates.
           Au final, on a gardé la logique de cette seconde approche parce qu'en XSLT, raisonner par templates et xsl:apply-templates colle vraiment à 
         la façon dont le langage est pensé dans le cours, sans empiler des conditions là où le filtrage se fait naturellement sur l'arbre, 
        et on a juste glissé normalize-space sur l'acte pour virer les retours à la ligne qui traînent dans actes.xml afin que la sortie reste
         propre et prête pour la suite (notamment la transformation vers le HTML du patient). -->
    <!--  Paramètre global : nom du patient (Alécole par défaut)    -->
    <xsl:param name="destinedName">Alécole</xsl:param>
    <!--  Accès aux actes NGAP dans actes.xml (même dossier que cabinet.xml)  -->
    <xsl:variable name="actes" select="document('actes.xml', /)/act:ngap"/>
    <!--  Template principal : point d'entrée sur la racine  -->
    <xsl:template match="/">
        <xsl:apply-templates select="cb:cabinet/cb:patients/cb:patient[cb:nom=$destinedName]"/>
    </xsl:template>
    <!--  Fiche du patient : état civil, adresse et visites triées par date  -->
    <xsl:template match="cb:patient">
        <patient>
            <nom>
                <xsl:value-of select="cb:nom"/>
            </nom>
            <prénom>
                <xsl:value-of select="cb:prénom"/>
            </prénom>
            <sexe>
                <xsl:value-of select="cb:sexe"/>
            </sexe>
            <naissance>
                <xsl:value-of select="cb:naissance"/>
            </naissance>
            <numéroSS>
                <xsl:value-of select="cb:numéro"/>
            </numéroSS>
            <xsl:apply-templates select="cb:adresse"/>
            <xsl:apply-templates select="cb:visite">
                <xsl:sort select="@date"/>
            </xsl:apply-templates>
        </patient>
    </xsl:template>
    <!--  Adresse : l'étage et le numéro ne sont écrits que s'ils existent  -->
    <xsl:template match="cb:adresse">
        <adresse>
            <xsl:apply-templates select="cb:étage"/>
            <xsl:apply-templates select="cb:numéro"/>
            <rue>
                <xsl:value-of select="cb:rue"/>
            </rue>
            <codePostal>
                <xsl:value-of select="cb:codePostal"/>
            </codePostal>
            <ville>
                <xsl:value-of select="cb:ville"/>
            </ville>
        </adresse>
    </xsl:template>
    <xsl:template match="cb:adresse/cb:étage">
        <étage>
            <xsl:value-of select="."/>
        </étage>
    </xsl:template>
    <xsl:template match="cb:adresse/cb:numéro">
        <numéro>
            <xsl:value-of select="."/>
        </numéro>
    </xsl:template>
    <!--  Une visite : sa date, son intervenant (s'il existe) et ses actes  -->
    <xsl:template match="cb:visite">
        <visite>
            <xsl:attribute name="date">
                <xsl:value-of select="@date"/>
            </xsl:attribute>
            <xsl:apply-templates select="@intervenant"/>
            <xsl:apply-templates select="cb:acte"/>
        </visite>
    </xsl:template>
    <!--  Intervenant : nom et prénom récupérés dans la liste des infirmiers  -->
    <xsl:template match="cb:visite/@intervenant">
        <xsl:variable name="id" select="."/>
        <xsl:variable name="infirmier" select="/cb:cabinet/cb:infirmiers/cb:infirmier[@id=$id]"/>
        <intervenant>
            <nom>
                <xsl:value-of select="$infirmier/cb:nom"/>
            </nom>
            <prénom>
                <xsl:value-of select="$infirmier/cb:prénom"/>
            </prénom>
        </intervenant>
    </xsl:template>
    <!--  Acte : libellé récupéré dans actes.xml via son identifiant  -->
    <xsl:template match="cb:acte">
        <xsl:variable name="id" select="@id"/>
        <acte>
            <xsl:value-of select="normalize-space($actes/act:actes/act:acte[@id=$id])"/>
        </acte>
    </xsl:template>
</xsl:stylesheet>