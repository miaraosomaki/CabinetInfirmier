using System.Xml;

namespace CabinetInfirmier.XML;

public static class CabinetXMLReader {

    //  on parcourt tout le document avec Read() et un switch sur le type de noeud

    static public void AnalyseGlobale(String filename) {
        XmlReader reader = XmlReader.Create(filename);
        // Read() ne renvoie jamais le noeud Document, on affiche donc le message avant la boucle
        Console.WriteLine("Entrée dans le document");
        while (reader.Read()) {
            switch (reader.NodeType) {
                case XmlNodeType.XmlDeclaration :
                    Console.WriteLine("Déclaration XML trouvée");
                    break;
                case XmlNodeType.Comment :
                    Console.WriteLine("Commentaire = <{0}>", reader.Value);
                    break;
                case XmlNodeType.Element :
                    Console.WriteLine("-> on entre dans l'élément {0} ({1} attributs)", reader.Name, reader.AttributeCount);
                    // on se déplace sur chaque attribut de l'élément, puis on remonte sur l'élément
                    for (int i = 0; i < reader.AttributeCount; i++) {
                        reader.MoveToAttribute(i);
                        Console.WriteLine("     -> un attribut {0} trouvé, de valeur {1}", reader.Name, reader.Value);
                    }
                    reader.MoveToElement();
                    // un élément vide (<acte ... />) n'a pas de balise de fin
                    if (reader.IsEmptyElement)
                        Console.WriteLine("<- on sort de l'élément {0}", reader.Name);
                    break;
                case XmlNodeType.Text :
                    Console.WriteLine("     du texte : {0}", reader.Value);
                    break;
                case XmlNodeType.EndElement :
                    Console.WriteLine("<- on sort de l'élément {0}", reader.Name);
                    break;
            } // end switch
        } // end while
        Console.WriteLine("Sortie du document");
    }

    // récupère le texte de toutes les balises qui s'appellent nomBalise
    // ex : GetTextes("./data/xml/cabinet.xml", "prénom") donne tous les prénoms
    static public List<String> GetTextes(String filename, String nomBalise) {
        XmlReader reader = XmlReader.Create(filename);
        List<String> textes = new List<String>();
        while (reader.Read()) {
            switch (reader.NodeType) {
                case XmlNodeType.Element :
                    if (reader.IsStartElement(nomBalise)) {
                        reader.Read(); // on passe sur le texte qui est dans la balise
                        textes.Add(reader.Value);
                    }
                    break;
            } // end switch
        } // end while
        return textes;
    }

    // pareil, mais seulement pour les balises nomBalise qui sont dans une balise nomParent
    // (il y a des <nom> partout : cabinet, infirmiers, patients)
    // ex : GetTextes("./data/xml/cabinet.xml", "nom", "infirmier") donne les noms des infirmiers
    static public List<String> GetTextes(String filename, String nomBalise, String nomParent) {
        XmlReader reader = XmlReader.Create(filename);
        List<String> textes = new List<String>();
        bool dansParent = false;
        while (reader.Read()) {
            switch (reader.NodeType) {
                case XmlNodeType.Element :
                    if (reader.Name == nomParent)
                        dansParent = true;
                    if (dansParent && reader.IsStartElement(nomBalise)) {
                        reader.Read();
                        textes.Add(reader.Value);
                    }
                    break;
                case XmlNodeType.EndElement :
                    if (reader.Name == nomParent)
                        dansParent = false;
                    break;
            } // end switch
        } // end while
        return textes;
    }

    // compte les actes différents (un HashSet évite les doublons), tous patients confondus
    static public int CountActesDifferents(String filename) {
        XmlReader reader = XmlReader.Create(filename);
        HashSet<String> ids = new HashSet<String>();
        while (reader.Read()) {
            switch (reader.NodeType) {
                case XmlNodeType.Element :
                    if (reader.IsStartElement("acte")) {
                        reader.MoveToFirstAttribute(); // le premier attribut de acte est id
                        ids.Add(reader.Value);
                    }
                    break;
            } // end switch
        } // end while
        return ids.Count;
    }

}